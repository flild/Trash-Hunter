using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    [Serializable]
    internal sealed class StoryFact
    {
        public string id;
        public int saveBit;
        public string textKey;
    }

    [Serializable]
    internal sealed class StoryCondition
    {
        public bool requiresSale;
        public string[] requiresFacts;
        public string[] excludesFacts;
        private int required;
        private int excluded;

        internal void Bind(StoryCatalog story)
        {
            required = story.Mask(requiresFacts);
            excluded = story.Mask(excludesFacts);
        }

        internal bool Allows(RunSnapshot run) => run != null &&
            (!requiresSale || run.hasSold) && (run.story & required) == required &&
            (excluded == 0 || (run.story & excluded) != excluded);
    }

    [Serializable]
    internal sealed class StoryEvidence
    {
        public string item;
        public bool secondYard;
        public string frontFact;
        public string backFact;
        public float inspectionPitch;
        public StoryCondition spawn;
        public string saleBlockKey;
        public string[] saleRequiresFacts;
        private int saleRequired;

        internal StoryFact Front { get; private set; }
        internal StoryFact Back { get; private set; }

        internal void Bind(StoryCatalog story)
        {
            Front = story.Fact(frontFact);
            Back = string.IsNullOrEmpty(backFact) ? null : story.Fact(backFact);
            spawn?.Bind(story);
            saleRequired = story.Mask(saleRequiresFacts);
        }

        internal StoryFact FactOn(bool reverse) => reverse ? Back : Front;

        internal bool CanSell(RunSnapshot run) =>
            saleRequired != 0 && (run.story & saleRequired) == saleRequired;
    }

    internal sealed class StoryCatalog
    {
        [Serializable]
        private sealed class Data
        {
            public StoryFact[] facts;
            public StoryEvidence[] evidence;
            public StoryCondition secondYard;
        }

        private readonly Dictionary<string, StoryFact> facts = new(StringComparer.Ordinal);
        private readonly Dictionary<string, StoryEvidence> evidence = new(StringComparer.Ordinal);
        private readonly StoryCondition secondYard;
        private readonly int knownBits;

        private StoryCatalog(Data data, LootCatalog loot)
        {
            foreach (var fact in data.facts)
            {
                if (string.IsNullOrWhiteSpace(fact?.id) || string.IsNullOrWhiteSpace(fact.textKey) ||
                    fact.saveBit <= 0 || (fact.saveBit & (fact.saveBit - 1)) != 0 ||
                    (knownBits & fact.saveBit) != 0 || !facts.TryAdd(fact.id, fact))
                    throw new InvalidOperationException("Invalid or duplicate story fact.");

                knownBits |= fact.saveBit;
            }

            foreach (var rule in data.evidence)
            {
                if (string.IsNullOrWhiteSpace(rule?.item) || !loot.OptionalLayoutKeys.Contains(rule.item) ||
                    string.IsNullOrWhiteSpace(rule.saleBlockKey) || !evidence.TryAdd(rule.item, rule))
                    throw new InvalidOperationException("Invalid or duplicate story evidence.");

                rule.Bind(this);
            }

            secondYard = data.secondYard;
            secondYard.Bind(this);
        }

        internal static StoryCatalog Load(LootCatalog loot) =>
            Parse(Resources.Load<TextAsset>("ChapterStory")?.text, loot);

        internal static StoryCatalog Parse(string json, LootCatalog loot)
        {
            var data = json == null ? null : JsonUtility.FromJson<Data>(json);
            if (data?.facts is not { Length: > 0 } || data.evidence == null || data.secondYard == null)
                throw new InvalidOperationException("ChapterStory is missing or invalid.");

            return new StoryCatalog(data, loot);
        }

        internal StoryFact Fact(string id)
        {
            if (id != null && facts.TryGetValue(id, out var fact))
                return fact;

            throw new InvalidOperationException($"Unknown story fact '{id}'.");
        }

        internal int Mask(string[] ids)
        {
            var mask = 0;
            if (ids != null)
                foreach (var id in ids)
                    mask |= Fact(id).saveBit;
            return mask;
        }

        internal StoryEvidence Evidence(string item) =>
            item != null && evidence.TryGetValue(item, out var rule) ? rule : null;

        internal bool CanVisitSecondYard(RunSnapshot run) => secondYard.Allows(run);

        internal string SaleBlock(RunSnapshot run, string item)
        {
            var rule = Evidence(item);
            return rule != null && !rule.CanSell(run) ? rule.saleBlockKey : null;
        }

        internal string ExpeditionEvidence(RunSnapshot run)
        {
            foreach (var rule in evidence.Values)
            {
                if (rule.secondYard == run.secondYard && rule.spawn?.Allows(run) != false &&
                    !Array.Exists(run.home, item => item.key == rule.item))
                    return rule.item;
            }

            return null;
        }

        internal bool ValidateSnapshot(RunSnapshot run)
        {
            // Authoring conditions apply to new actions. Published facts and visits
            // remain valid after a requirement changes.
            return (run.story & ~knownBits) == 0 &&
                (!run.secondYard || (run.location == RunLocation.Search && run.pileGeneratorVersion >= 3)) &&
                !Array.Exists(run.world, item => Evidence(item.key) is { } rule && rule.secondYard != run.secondYard);
        }
    }
}
