using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace TrashHunter
{
    internal static class PileSelection
    {
        private sealed class Candidate
        {
            internal LootCatalog.Entry Entry;
            internal int Group, Form, Condition, Weight;
            internal string[] Brands;
            internal Vector3 Size;
        }

        // Two saleable singles at the front, then the contents of the shells, then loose stock.
        internal static List<WorldItem> Draw(PileRules rules, PileRules.Stage stage, int grade,
            IEnumerable<SearchItem> items, Random random, int pileVersion = int.MaxValue)
        {
            var profile = stage.settings;
            var batch = profile.batches[grade];
            var tiers = (int[])batch.tiers.Clone();
            var forms = (int[])batch.forms.Clone();
            var condition = (int[])batch.condition.Clone();
            var weights = (stage.modelWeights ?? Array.Empty<PileRules.Weight>()).ToDictionary(w => w.model, w => w.weight);
            var pool = new List<Candidate>();
            foreach (var item in items.OrderBy(view => view.Id, StringComparer.Ordinal))
            {
                var entry = item.Entry;
                if (item.OptionalLayout || item.LegacyLayoutOnly || item.IsPackage || ItemCache.IsFind(item.Id) ||
                    entry.introducedInPile > pileVersion || entry.Definition.Price <= 0) continue;
                var group = rules.Category(entry.modelId);
                if (group < 0 || profile.categories[group] == 0) continue;
                var weight = weights.TryGetValue(entry.modelId, out var custom) ? custom : 1;
                if (weight == 0) continue;
                var cells = entry.size.x * entry.size.y;
                pool.Add(new Candidate
                {
                    Entry = entry, Form = cells <= 2 ? 0 : cells <= 6 ? 1 : 2, Group = group, Weight = weight,
                    Condition = rules.Condition(entry), Brands = entry.Brands().ToArray(),
                    Size = item.GetComponent<BoxCollider>().size
                });
            }

            var count = forms.Sum();
            var result = new List<WorldItem>(count);
            var models = new HashSet<string>();
            var washable = new List<int>();
            for (int index = 0; index < count; index++)
            {
                var package = index is 2 or 3 ? "sack-a" : index == 4 && profile.parcel ? "parcel-a" : null;
                var reserve = index < 2;
                var restricted = reserve || package != null;
                // Resolve scarce large and medium shapes before filling the remaining small positions.
                var form = restricted ? 0 : Array.FindLastIndex(forms, n => n > 0);
                var eligible = pool.Where(c => (!reserve || c.Entry.size == Vector2Int.one) &&
                    (package == null || Fits(c, package)) &&
                    (models.Count + count - index > profile.minimumModels || !models.Contains(c.Entry.modelId))).ToList();
                if (eligible.Count == 0) throw new InvalidDataException($"PileGeneration: {stage.id}, position {index}");
                if (!restricted && !eligible.Any(c => c.Form == form))
                    form = eligible.OrderBy(c => Math.Abs(c.Form - form)).First().Form;
                if (!restricted) eligible.RemoveAll(c => c.Form != form);

                var options = new List<(Candidate Item, string Brand, int Tier, double Score)>();
                var counts = new int[profile.categories.Length];
                foreach (var candidate in eligible)
                {
                    var entry = candidate.Entry;
                    counts[candidate.Group]++;
                    foreach (var brand in candidate.Brands)
                    {
                        var tier = entry.TierFor(brand);
                        var value = entry.BaseValueFor(brand) - entry.conditionDiscount;
                        if (reserve && value <= entry.heavyDirtDiscount) continue;
                        double score = candidate.Weight * (condition[candidate.Condition] > 0 ? 5 : 1);
                        score *= tiers[tier - 1] > 0 ? 40 : 1;
                        if (tiers[4] > 0 && tier == 4) score *= 2;
                        if (models.Contains(entry.modelId)) score *= .12;
                        if (entry.heavyDirtDiscount > 0 && washable.Count < batch.dirt[2]) score *= 2;
                        score /= candidate.Brands.Length;
                        options.Add((candidate, brand, tier, score));
                    }
                }
                if (options.Count == 0) throw new InvalidDataException($"PileGeneration: no saleable item in {stage.id}");
                // Category mass is independent of the number of models and brand variants in the group.
                double Weight(int group, double score) => score * profile.categories[group] / counts[group];
                var roll = random.NextDouble() * options.Sum(o => Weight(o.Item.Group, o.Score));
                var chosen = options.First(o => (roll -= Weight(o.Item.Group, o.Score)) <= 0);
                var selected = chosen.Item;
                pool.Remove(selected);
                models.Add(selected.Entry.modelId);
                forms[restricted ? 0 : Array.FindLastIndex(forms, n => n > 0)]--;
                condition[selected.Condition]--;
                tiers[chosen.Tier - 1]--;
                if (selected.Entry.heavyDirtDiscount > 0) washable.Add(index);
                result.Add(new WorldItem { key = selected.Entry.id, brandId = chosen.Brand,
                    package = package, originalPackage = package });
            }

            // Non-washable models are always clean. Sample without replacement among the rest.
            var heavy = batch.dirt[2];
            var light = batch.dirt[1];
            foreach (var index in washable.OrderBy(_ => random.Next()))
            {
                var item = result[index];
                item.dirt = heavy-- > 0 ? DirtLevel.Heavy : light-- > 0 ? DirtLevel.Light : DirtLevel.Clean;
                result[index] = item;
            }
            return result;
        }

        private static bool Fits(Candidate candidate, string shell)
        {
            if (candidate.Form != 0) return false;
            var size = candidate.Size;
            // Two separate layers inside the sack, one inside the rigid box.
            if (shell == "sack-a")
                return candidate.Group == 0 && size.x <= .44f && size.z <= .35f && size.y <= .15f;
            return size.x <= .51f && size.z <= .37f && size.y <= .25f;
        }
    }
}
