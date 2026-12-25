using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace TrashHunter
{
    // Order in the file is significant: the last unlocked stage wins.
    [Serializable]
    internal sealed class PileRules
    {
        [Serializable] internal sealed class Stage
        {
            public string id, profile;
            public int fromExpedition;
            public bool requiresSale;
            public string[] requiresFacts;
            public int[] chances;
            public Weight[] modelWeights = Array.Empty<Weight>();
            [NonSerialized] internal int facts;
            [NonSerialized] internal Profile settings;
        }

        [Serializable] internal sealed class Weight { public string model; public int weight; }
        [Serializable] internal sealed class Group { public string[] models; }
        [Serializable] internal sealed class Profile
        {
            public string id;
            public bool parcel;
            public int minimumModels;
            public int[] categories;
            public Batch[] batches;
        }

        [Serializable] internal sealed class Batch
        {
            public int[] tiers, forms, condition, dirt;
        }

        [Serializable] internal sealed class EventRule
        {
            public string id, smallProfile, largeProfile;
            public int weight;
            [NonSerialized] internal ExpeditionEvent kind;
            [NonSerialized] internal Profile small, large;
        }

        public Stage[] stages;
        public Profile[] profiles;
        public Group[] groups;
        public string[] damaged, worn;
        public int ordinaryEventWeight, leadChancePercent;
        public EventRule[] events;

        internal static PileRules Load(StoryCatalog story, LootCatalog catalog) =>
            Parse(Resources.Load<TextAsset>("PileGeneration")?.text, story, catalog);

        internal static PileRules Parse(string json, StoryCatalog story, LootCatalog catalog)
        {
            var rules = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<PileRules>(json);
            if (rules?.stages is not { Length: > 0 } || rules.profiles is not { Length: > 0 } ||
                rules.groups is not { Length: > 0 } || rules.damaged == null || rules.worn == null)
                throw Invalid("root");

            var models = new HashSet<string>();
            var available = catalog.LayoutKeys.Select(key => catalog[key].modelId).ToHashSet();
            foreach (var group in rules.groups)
            {
                if (group?.models == null || group.models.Any(id => !available.Contains(id) || !models.Add(id)))
                    throw Invalid("groups");
            }
            if (rules.damaged.Concat(rules.worn).Any(id => !catalog.LayoutKeys.Contains(id)) ||
                rules.damaged.Intersect(rules.worn).Any()) throw Invalid("condition");

            var profiles = new Dictionary<string, Profile>();
            foreach (var profile in rules.profiles)
            {
                if (profile == null || string.IsNullOrWhiteSpace(profile.id) || !profiles.TryAdd(profile.id, profile) ||
                    !Valid(profile.categories, rules.groups.Length) || profile.batches is not { Length: 3 })
                    throw Invalid("profiles");
                foreach (var batch in profile.batches)
                {
                    if (batch == null || !Valid(batch.tiers, 5) || !Valid(batch.forms, 3) ||
                        !Valid(batch.condition, 3) || !Valid(batch.dirt, 3)) throw Invalid(profile.id);
                    var count = batch.forms.Sum();
                    if (count < (profile.parcel ? 5 : 4) || count > 16 || batch.forms[0] < (profile.parcel ? 5 : 4) ||
                        profile.minimumModels < 1 || profile.minimumModels > count ||
                        batch.tiers.Sum() != count || batch.condition.Sum() != count || batch.dirt.Sum() != count)
                        throw Invalid(profile.id);
                }
            }

            var ids = new HashSet<string>();
            foreach (var stage in rules.stages)
            {
                if (stage == null || string.IsNullOrWhiteSpace(stage.id) || !ids.Add(stage.id) ||
                    string.IsNullOrEmpty(stage.profile) || !profiles.TryGetValue(stage.profile, out stage.settings) ||
                    stage.fromExpedition < 0 || !Valid(stage.chances, 3)) throw Invalid("stages");
                if (stage.requiresFacts != null && stage.requiresFacts.Any(string.IsNullOrEmpty))
                    throw Invalid(stage.id);
                stage.facts = story.Mask(stage.requiresFacts);
                var weighted = new HashSet<string>();
                foreach (var weight in stage.modelWeights ?? Array.Empty<Weight>())
                    if (weight == null || !models.Contains(weight.model) || !weighted.Add(weight.model) ||
                        weight.weight is < 0 or > 1000) throw Invalid(stage.id);
            }
            var initial = rules.stages[0];
            if (initial.fromExpedition > 1 || initial.facts != 0 || initial.requiresSale) throw Invalid(initial.id);
            if (rules.ordinaryEventWeight is < 1 or > 10000 || rules.leadChancePercent is < 0 or > 100 ||
                rules.events == null || rules.events.Length != Enum.GetValues(typeof(ExpeditionEvent)).Length - 1)
                throw Invalid("events");
            var eventIds = new HashSet<ExpeditionEvent>();
            foreach (var item in rules.events)
            {
                if (item == null || !Enum.TryParse(item.id, out item.kind) || item.kind == ExpeditionEvent.None ||
                    !Enum.IsDefined(typeof(ExpeditionEvent), item.kind) || !eventIds.Add(item.kind) ||
                    item.weight is < 0 or > 10000 || string.IsNullOrEmpty(item.smallProfile) ||
                    string.IsNullOrEmpty(item.largeProfile) || !profiles.TryGetValue(item.smallProfile, out item.small) ||
                    !profiles.TryGetValue(item.largeProfile, out item.large)) throw Invalid("events");
            }
            return rules;
        }

        private static bool Valid(int[] values, int count) => values?.Length == count &&
            values.All(value => value is >= 0 and <= 10000) && values.Any(value => value > 0);

        private static InvalidDataException Invalid(string field) => new($"PileGeneration.json: {field}");

        internal Stage Resolve(RunSnapshot run)
        {
            var stage = stages.Last(candidate => run.expedition >= candidate.fromExpedition &&
                (!candidate.requiresSale || run.hasSold) && (run.story & candidate.facts) == candidate.facts);
            if (run.pileEvent == ExpeditionEvent.None) return stage;
            var selected = events.Single(item => item.kind == run.pileEvent);
            return new Stage { id = stage.id, chances = stage.chances, modelWeights = stage.modelWeights,
                settings = stage.settings.parcel ? selected.large : selected.small };
        }

        internal static bool AllowsEvent(int expedition, SearchYard yard) =>
            expedition >= 5 && yard != SearchYard.Starter;

        internal ExpeditionEvent RollEvent(int seed, int expedition, SearchYard yard)
        {
            if (!AllowsEvent(expedition, yard)) return ExpeditionEvent.None;
            var random = new Random(unchecked(seed ^ (0x4D2B7931 + (int)yard * 104729)));
            var roll = random.Next(ordinaryEventWeight + events.Sum(item => item.weight));
            if (roll < ordinaryEventWeight) return ExpeditionEvent.None;
            roll -= ordinaryEventWeight;
            foreach (var item in events)
                if ((roll -= item.weight) < 0) return item.kind;
            throw Invalid("events");
        }

        internal int Condition(LootCatalog.Entry entry) => damaged.Contains(entry.id) ? 2 :
            entry.conditionDiscount != 0 || worn.Contains(entry.id) ? 1 : 0;

        internal int Category(string model) => Array.FindIndex(groups, group => group.models.Contains(model));

        internal static int Roll(Random random, int[] weights)
        {
            var roll = random.Next(weights.Sum());
            for (int i = 0; i < weights.Length; i++)
                if ((roll -= weights[i]) < 0) return i;
            throw Invalid("weights");
        }
    }
}
