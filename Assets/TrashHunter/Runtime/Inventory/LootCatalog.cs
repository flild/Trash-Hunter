using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    internal enum BenchCheck { None, Working, LampHinge, Specialist, RadioDial, LampPower }

    internal sealed class LootCatalog
    {
        [Serializable]
        internal sealed class Entry
        {
            public string id;
            public string name;
            public int tier;
            public string modelId;
            public SprayColor sprayColor;
            public string brandId;
            public bool fixedBrand;
            public bool brandMarkingUnreadable;
            public int conditionDiscount;
            public int lightDirtDiscount;
            public int heavyDirtDiscount;
            public BenchCheck benchCheck;
            public string repairPart;
            public string salvagePart;
            public int scrapValue;
            public int specialistFee;
            public int specialistSaleValue;
            public string specialistCondition;
            public string condition;
            public int introducedInStoryPile;
            public Vector2Int size;
            public string[] packingShape;
            public Vector3 packingEuler;
            public Vector3 inspectionEuler;
            public bool legacyLayoutOnly;
            public bool optionalLayout;
            public bool firstYardOnly;
            public int introducedInPile;
            public string[] contents = Array.Empty<string>();

            private Model model;
            private BagFootprint? packingFootprint;

            public string DefaultBrandId => string.IsNullOrEmpty(brandId) ? model.ReferenceBrandId : brandId;
            public string ModelCode => model.code;
            public int ReferenceValue => model.baseValue;
            public LootDefinition Definition => new(name, tier, ReferenceValue, conditionDiscount, condition, size, packingFootprint);

            internal void Bind(Model sharedModel)
            {
                model = sharedModel;
                if (packingShape != null)
                {
                    if (size.x <= 0 || size.y <= 0)
                        throw new InvalidOperationException($"Loot '{id}' cannot have a packing shape without a carry size.");
                    try
                    {
                        packingFootprint = new BagFootprint(packingShape);
                    }
                    catch (ArgumentException exception)
                    {
                        throw new InvalidOperationException($"Invalid packing shape on loot '{id}'.", exception);
                    }
                }
                if (!AcceptsBrand(DefaultBrandId) || fixedBrand && string.IsNullOrEmpty(DefaultBrandId))
                    throw new InvalidOperationException($"Invalid default brand on loot '{id}'.");
                if (specialistSaleValue < 0 || specialistSaleValue > ReferenceValue)
                    throw new InvalidOperationException($"Invalid specialist sale value on loot '{id}'.");
                if (scrapValue < 0 || scrapValue > ReferenceValue || (scrapValue > 0) != !string.IsNullOrEmpty(salvagePart))
                    throw new InvalidOperationException($"Invalid salvage data on loot '{id}'.");
            }

            public bool AcceptsBrand(string assignedBrandId) => model.AcceptsBrand(assignedBrandId) &&
                (!fixedBrand || assignedBrandId == DefaultBrandId);

            internal IEnumerable<string> Brands()
            {
                yield return DefaultBrandId;
                if (fixedBrand) yield break;
                if (model.ReferenceBrandId != DefaultBrandId) yield return model.ReferenceBrandId;
                foreach (var alternate in model.alternateBrandIds)
                    if (alternate != DefaultBrandId) yield return alternate;
            }

            public Brand BrandFor(string assignedBrandId) => model.BrandFor(assignedBrandId);

            public int TierFor(string assignedBrandId) => BrandFor(assignedBrandId)?.tier ?? model.UnbrandedTier;

            public int BaseValueFor(string assignedBrandId) => model.BaseValueFor(assignedBrandId);

            public int DirtDiscount(DirtLevel dirt) => dirt switch
            {
                DirtLevel.Light => lightDirtDiscount,
                DirtLevel.Heavy => heavyDirtDiscount,
                _ => 0
            };
        }

        [Serializable]
        internal sealed class Brand
        {
            public string id;
            public string nameRu;
            public string nameEn;
            public string mark;
            public int tier;
        }

        [Serializable]
        internal sealed class Model
        {
            public string id;
            public string code;
            public int baseValue;
            public bool outsideTiers;
            public string referenceBrandId;
            public string[] alternateBrandIds = Array.Empty<string>();

            private readonly Dictionary<string, (Brand Brand, int BaseValue)> variants = new(StringComparer.Ordinal);

            public string ReferenceBrandId => string.IsNullOrEmpty(referenceBrandId) ? null : referenceBrandId;
            public int UnbrandedTier => outsideTiers ? 0 : 1;

            public void Bind(IReadOnlyDictionary<string, Brand> brands, int[] percentages)
            {
                if (baseValue < 0 || alternateBrandIds == null)
                    throw new InvalidOperationException($"Invalid data for loot model '{id}'.");
                if (ReferenceBrandId == null)
                {
                    if (alternateBrandIds.Length > 0)
                        throw new InvalidOperationException($"Loot model '{id}' needs a reference brand.");
                    return;
                }

                if (outsideTiers || baseValue == 0 || !brands.TryGetValue(ReferenceBrandId, out var reference))
                    throw new InvalidOperationException($"Invalid reference brand on loot model '{id}'.");

                variants.Add(reference.id, (reference, baseValue));
                foreach (var brandId in alternateBrandIds)
                {
                    if (string.IsNullOrEmpty(brandId) || !brands.TryGetValue(brandId, out var brand) ||
                        variants.ContainsKey(brandId))
                        throw new InvalidOperationException($"Invalid alternate brand '{brandId}' on loot model '{id}'.");

                    var scaled = (decimal)baseValue * percentages[brand.tier - 2] / percentages[reference.tier - 2];
                    var value = 10 * (int)Math.Round(scaled / 10, MidpointRounding.AwayFromZero);
                    variants.Add(brandId, (brand, value));
                }
            }

            public bool AcceptsBrand(string brandId) => string.IsNullOrEmpty(brandId)
                ? ReferenceBrandId == null
                : variants.ContainsKey(brandId);

            public Brand BrandFor(string brandId) => string.IsNullOrEmpty(brandId) ? null : variants[brandId].Brand;

            public int BaseValueFor(string brandId) => string.IsNullOrEmpty(brandId) ? baseValue : variants[brandId].BaseValue;
        }

        [Serializable]
        private sealed class Data
        {
            public int[] brandTierPercentages = Array.Empty<int>();
            public Brand[] brands = Array.Empty<Brand>();
            public Model[] models = Array.Empty<Model>();
            public Entry[] items = Array.Empty<Entry>();
        }

        private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);

        public HashSet<string> LayoutKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> SecondYardKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> OptionalLayoutKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> PackageKeys { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> InitialPackages { get; } = new(StringComparer.Ordinal);

        private LootCatalog(Data data)
        {
            var percentages = data.brandTierPercentages;
            if (percentages is not { Length: 4 } || percentages[0] <= 0 ||
                percentages[0] >= percentages[1] || percentages[1] >= percentages[2] || percentages[2] >= percentages[3])
                throw new InvalidOperationException("LootCatalog needs increasing percentages for brand tiers 2 through 5.");

            var brands = new Dictionary<string, Brand>(StringComparer.Ordinal);
            foreach (var brand in data.brands)
            {
                if (brand == null || string.IsNullOrWhiteSpace(brand.id) || brand.tier is < 2 or > 5 ||
                    string.IsNullOrWhiteSpace(brand.nameRu) || string.IsNullOrWhiteSpace(brand.nameEn) ||
                    string.IsNullOrWhiteSpace(brand.mark) || !brands.TryAdd(brand.id, brand))
                    throw new InvalidOperationException($"Invalid or duplicate loot brand '{brand?.id}'.");
            }

            var models = new Dictionary<string, Model>(StringComparer.Ordinal);
            foreach (var model in data.models)
            {
                if (model == null || string.IsNullOrWhiteSpace(model.id) || !models.TryAdd(model.id, model))
                    throw new InvalidOperationException($"Invalid or duplicate loot model '{model?.id}'.");
                model.Bind(brands, percentages);
            }

            foreach (var item in data.items)
            {
                if (item == null || string.IsNullOrEmpty(item.modelId) || !models.TryGetValue(item.modelId, out var model))
                    throw new InvalidOperationException($"Invalid model on loot '{item?.id}'.");
                item.Bind(model);
                entries.Add(item.id, item);
                if (item.contents.Length > 0)
                {
                    PackageKeys.Add(item.id);
                    foreach (var id in item.contents)
                        InitialPackages.Add(id, item.id);
                }
                else if (item.optionalLayout)
                    OptionalLayoutKeys.Add(item.id);
                else if (!item.legacyLayoutOnly && !ItemCache.IsFind(item.id))
                {
                    LayoutKeys.Add(item.id);
                    if (!item.firstYardOnly)
                        SecondYardKeys.Add(item.id);
                }
            }

            foreach (var id in InitialPackages.Keys)
                if (!SecondYardKeys.Contains(id))
                    throw new InvalidOperationException($"Invalid package content in LootCatalog: '{id}'.");
            foreach (var item in entries.Values)
                if (!string.IsNullOrEmpty(item.salvagePart) &&
                    (!entries.ContainsKey(item.salvagePart) || !IsWorkbenchPart(item.salvagePart)))
                    throw new InvalidOperationException($"Invalid salvage part on loot '{item.id}'.");
        }

        public static LootCatalog Load() => Parse(Resources.Load<TextAsset>("LootCatalog")?.text);

        internal static LootCatalog Parse(string json)
        {
            var data = json != null ? JsonUtility.FromJson<Data>(json) : null;
            if (data?.items is not { Length: > 0 } || data.models is not { Length: > 0 } ||
                data.brands == null)
                throw new InvalidOperationException("LootCatalog is missing or empty.");

            return new LootCatalog(data);
        }

        public Entry this[string id] => entries[id];

        internal IEnumerable<string> FirstYardKeys(int pileVersion) =>
            LayoutKeys.Where(id => entries[id].introducedInPile <= pileVersion);

        internal string DefaultBrandFor(string id) =>
            !string.IsNullOrEmpty(id) && entries.TryGetValue(id, out var item) ? item.DefaultBrandId : null;

        internal static bool IsRadioDial(string id) => id is "dial-a" or "dial-b";
        internal static bool IsWorkbenchPart(string id) => IsRadioDial(id) || id is "strip-a" or "strip-b" or "plug-a" or "plug-b";

        public bool TryGetDefinition(string id, out LootDefinition definition)
        {
            var found = entries.TryGetValue(id, out var item);
            definition = found ? item.Definition : default;
            return found;
        }
    }
}
