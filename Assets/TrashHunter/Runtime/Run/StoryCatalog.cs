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
    internal sealed class StoryJournalGoal
    {
        public string textKey;
        public StoryCondition condition;
    }

    [Serializable]
    internal sealed class StoryEvidence
    {
        public string item;
        public bool secondYard;
        public string frontFact;
        public string backFact;
        public string recordingFact;
        public float inspectionPitch;
        public StoryCondition spawn;
        public string saleBlockKey;
        public string[] saleRequiresFacts;
        private int saleRequired;

        internal StoryFact Front { get; private set; }
        internal StoryFact Back { get; private set; }
        internal StoryFact Recording { get; private set; }

        internal void Bind(StoryCatalog story)
        {
            Front = story.Fact(frontFact);
            Back = string.IsNullOrEmpty(backFact) ? null : story.Fact(backFact);
            Recording = string.IsNullOrEmpty(recordingFact) ? null : story.Fact(recordingFact);
            if (Recording != null && (Recording == Front || Recording == Back))
                throw new InvalidOperationException("The recording must grant a different fact from the visible sides.");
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
            public StoryJournalGoal[] journalGoals;
        }

        private readonly Dictionary<string, StoryFact> facts = new(StringComparer.Ordinal);
        private readonly Dictionary<string, StoryEvidence> evidence = new(StringComparer.Ordinal);
        private readonly StoryFact[] factsInOrder;
        private readonly StoryEvidence[] evidenceInOrder;
        private readonly StoryJournalGoal[] journalGoals;
        private readonly StoryCondition secondYard;
        private readonly int knownBits;

        private StoryCatalog(Data data, LootCatalog loot)
        {
            factsInOrder = data.facts;
            evidenceInOrder = data.evidence;
            for (var i = 0; i < data.facts.Length; i++)
            {
                var fact = data.facts[i];
                if (string.IsNullOrWhiteSpace(fact?.id) || string.IsNullOrWhiteSpace(fact.textKey))
                    throw new InvalidOperationException($"facts[{i}] ('{fact?.id}'): missing ID or text key.");
                if (facts.ContainsKey(fact.id))
                    throw new InvalidOperationException($"facts[{i}] ('{fact.id}'): duplicate ID.");
                if (fact.saveBit <= 0 || (fact.saveBit & (fact.saveBit - 1)) != 0 || (knownBits & fact.saveBit) != 0)
                    throw new InvalidOperationException($"facts[{i}] ('{fact.id}'): invalid or occupied saveBit {fact.saveBit}.");

                facts.Add(fact.id, fact);
                knownBits |= fact.saveBit;
            }

            for (var i = 0; i < data.evidence.Length; i++)
            {
                var rule = data.evidence[i];
                if (string.IsNullOrWhiteSpace(rule?.item) || !loot.OptionalLayoutKeys.Contains(rule.item) ||
                    string.IsNullOrWhiteSpace(rule.saleBlockKey))
                    throw new InvalidOperationException($"evidence[{i}] ('{rule?.item}'): invalid item or sale text key.");
                if (!evidence.TryAdd(rule.item, rule))
                    throw new InvalidOperationException($"evidence[{i}] ('{rule.item}'): duplicate item ID.");

                try
                {
                    rule.Bind(this);
                    if (rule.Recording != null && loot[rule.item].specialistFee <= 0)
                        throw new InvalidOperationException("The recording requires an available specialist repair.");
                }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException($"evidence[{i}] ('{rule.item}'): {error.Message}", error);
                }
            }

            secondYard = data.secondYard;
            try
            {
                secondYard.Bind(this);
            }
            catch (InvalidOperationException error)
            {
                throw new InvalidOperationException($"secondYard: {error.Message}", error);
            }

            journalGoals = data.journalGoals ?? Array.Empty<StoryJournalGoal>();
            for (var i = 0; i < journalGoals.Length; i++)
            {
                var goal = journalGoals[i];
                if (goal?.condition == null || goal.textKey == null ||
                    (goal.textKey.Length > 0 && string.IsNullOrWhiteSpace(goal.textKey)))
                    throw new InvalidOperationException($"journalGoals[{i}]: missing condition or invalid text key.");

                try
                {
                    goal.condition.Bind(this);
                }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException($"journalGoals[{i}]: {error.Message}", error);
                }
            }
        }

        internal static StoryCatalog Load(LootCatalog loot) =>
            Parse(Resources.Load<TextAsset>("ChapterStory")?.text, loot);

        internal static StoryCatalog Parse(string json, LootCatalog loot)
        {
            var data = json == null ? null : JsonUtility.FromJson<Data>(json);
            if (data?.facts is not { Length: > 0 })
                throw new InvalidOperationException("facts: missing fact definitions.");
            if (data.evidence == null)
                throw new InvalidOperationException("evidence: missing evidence list.");
            if (data.secondYard == null)
                throw new InvalidOperationException("secondYard: missing yard transition.");

            return new StoryCatalog(data, loot);
        }

        internal IEnumerable<StoryFact> Facts => factsInOrder;
        internal IEnumerable<StoryEvidence> EvidenceRules => evidenceInOrder;
        internal IReadOnlyList<StoryJournalGoal> JournalGoals => journalGoals;

        internal string JournalGoal(RunSnapshot run)
        {
            foreach (var goal in journalGoals)
                if (goal.condition.Allows(run))
                    return goal.textKey.Length == 0 ? null : goal.textKey;

            return null;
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
            if (run.residentialYard || run.starterYard)
                return null;
            // One place per visit. Chapter order gives new leads priority over repeat finds.
            foreach (var rule in evidenceInOrder)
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
                !Array.Exists(run.world, item => Evidence(item.key) is { } rule &&
                    (run.residentialYard || run.starterYard || rule.secondYard != run.secondYard));
        }
    }
}
