using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace TrashHunter.Authoring
{
    public static class StoryEpisodeDiagnostics
    {
        private const string StoryFile = "ChapterStory.json";
        private const string DialogueFile = "TraderDialogue.json";

        // Published fact bits are stored in autosaves.
        private static readonly (string Id, int Bit)[] PublishedFacts =
        {
            ("house-address", 1),
            ("tag-batch", 2),
            ("workshop-lead", 4),
            ("recorder-batch", 8),
            ("recorder-recording", 16),
            ("recycling-plant", 32),
            ("childhood-friend", 64)
        };

        public static string Check() => Check(StoryEpisodeDocument.ResourceFolder);

        public static string Check(string resourceFolder)
        {
            var folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), resourceFolder);
            var loot = ReadCatalog(folder, "LootCatalog.json", (json, _) => LootCatalog.Parse(json));
            var story = ReadCatalog(folder, StoryFile, (json, document) =>
            {
                // JsonUtility can supply an empty condition when this property is omitted.
                if (document["secondYard"] is not JObject)
                    throw new InvalidOperationException("secondYard: отсутствует условие перехода во двор.");
                if (document["journalGoals"] is JArray goals)
                    for (var i = 0; i < goals.Count; i++)
                        if (goals[i] is not JObject goal || goal["condition"] is not JObject ||
                            goal["textKey"]?.Type != JTokenType.String)
                            throw new InvalidOperationException($"journalGoals[{i}]: проверьте condition и textKey.");

                return StoryCatalog.Parse(json, loot);
            });
            var quests = ReadCatalog(folder, "QuestCatalog.json", (json, _) => QuestCatalog.Parse(json, loot));
            var dialogue = ReadCatalog(folder, DialogueFile, (json, _) => DialogueCatalog.Parse(json, quests, story));

            var errors = new List<string>();
            var facts = story.Facts.ToDictionary(fact => fact.id, StringComparer.Ordinal);
            var evidence = story.EvidenceRules.ToArray();
            foreach (var (id, bit) in PublishedFacts)
                if (!facts.TryGetValue(id, out var fact) || fact.saveBit != bit)
                    errors.Add(Message(StoryFile, $"facts['{id}']: автослоты требуют saveBit {bit}."));

            CheckTextKeys(folder, story, evidence, dialogue.Topics, errors);
            CheckReachability(story, quests, dialogue.Topics, evidence, errors);

            if (errors.Count > 0)
                throw new InvalidOperationException(string.Join(Environment.NewLine, errors));

            return $"Глава 1: проверены факты ({facts.Count}), вещдоки ({evidence.Length}), темы " +
                $"({dialogue.Topics.Count}) и переход secondYard.";
        }

        private static T ReadCatalog<T>(string folder, string file, Func<string, JObject, T> parse)
        {
            try
            {
                var json = File.ReadAllText(Path.Combine(folder, file));
                var document = JObject.Parse(json,
                    new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                return parse(json, document);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or
                JsonException or ArgumentException or InvalidOperationException)
            {
                throw new InvalidOperationException(Message(file, error.Message), error);
            }
        }

        private static string Message(string file, string detail) => $"Глава 1 · {file} · {detail}";

        private static void CheckTextKeys(string folder, StoryCatalog story,
            StoryEvidence[] evidence, IReadOnlyList<DialogueTopic> topics, List<string> errors)
        {
            foreach (var locale in new[] { "ru", "en" })
            {
                var file = $"Localization/{locale}.json";
                var keys = ReadCatalog(folder, file, (_, document) =>
                {
                    if (document["entries"] is not JArray entries)
                        throw new InvalidOperationException("entries: отсутствует список строк.");

                    return entries.OfType<JObject>()
                        .Where(entry => !string.IsNullOrWhiteSpace(entry.Value<string>("value")))
                        .Values<string>("key").ToHashSet(StringComparer.Ordinal);
                });

                foreach (var fact in story.Facts)
                    CheckKey(StoryFile, $"facts['{fact.id}'].textKey", fact.textKey);
                for (var i = 0; i < story.JournalGoals.Count; i++)
                {
                    var key = story.JournalGoals[i].textKey;
                    if (key.Length > 0)
                        CheckKey(StoryFile, $"journalGoals[{i}].textKey", key);
                }
                foreach (var rule in evidence)
                    CheckKey(StoryFile, $"evidence['{rule.item}'].saleBlockKey", rule.saleBlockKey);
                foreach (var topic in topics)
                {
                    var record = $"topics['{topic.id}']";
                    CheckKey(DialogueFile, record + ".textKey", topic.textKey);
                    CheckKey(DialogueFile, record + ".replyKey", topic.replyKey);
                    if (topic.action == DialogueAction.RecordStoryFact)
                    {
                        CheckKey(DialogueFile, record + ".confirmKey", topic.confirmKey);
                        CheckKey(DialogueFile, record + ".failureKey", topic.failureKey);
                    }
                }

                void CheckKey(string catalog, string field, string key)
                {
                    if (!keys.Contains(key))
                        errors.Add(Message(catalog, $"{field}: ключ '{key}' отсутствует в {file}."));
                }
            }
        }

        private static void CheckReachability(StoryCatalog story, QuestCatalog quests,
            IReadOnlyList<DialogueTopic> topics, StoryEvidence[] evidence, List<string> errors)
        {
            var pendingTopics = topics.Select(topic => topic.id).ToHashSet(StringComparer.Ordinal);
            var pendingEvidence = evidence.Select(rule => rule.item).ToHashSet(StringComparer.Ordinal);
            var producedFacts = evidence.SelectMany(rule => new[] { rule.Front, rule.Back, rule.Recording })
                .Concat(topics.Select(topic => topic.GrantedFact)).Where(fact => fact != null)
                .Aggregate(0, (mask, fact) => mask | fact.saveBit);
            var evidenceBits = evidence.Select((rule, i) => (rule.item, Bit: BigInteger.One << i))
                .ToDictionary(entry => entry.item, entry => entry.Bit, StringComparer.Ordinal);
            var pendingFacts = producedFacts;
            var secondYardReached = false;

            // Each queued state is one attainable combination. Merging facts from
            // different paths would give wrong answers for excludesFacts.
            var queue = new Queue<(int Facts, bool Sold, BigInteger Stock)>();
            var visited = new HashSet<(int Facts, bool Sold, BigInteger Stock)>();
            Enqueue(0, false, BigInteger.Zero);
            while (queue.TryDequeue(out var state))
            {
                pendingFacts &= ~state.Facts;
                var run = new RunSnapshot { story = state.Facts, hasSold = state.Sold };
                // The first yard supplies ordinary loot that can be sold before any story step.
                if (!state.Sold)
                    Enqueue(state.Facts, true, state.Stock);

                foreach (var topic in topics)
                {
                    // Accepting an optional quest cannot unlock facts. Reachability
                    // considers the branch where its offer is still available.
                    if ((!string.IsNullOrEmpty(topic.availableQuestId) &&
                        quests.TryGet(topic.availableQuestId, out var quest) && quest.requiresSale && !state.Sold) ||
                        topic.condition?.Allows(run) == false)
                        continue;

                    var fact = topic.GrantedFact;
                    if (fact != null && (state.Facts & fact.saveBit) != 0)
                        continue;

                    pendingTopics.Remove(topic.id);
                    if (fact != null)
                        Enqueue(state.Facts | fact.saveBit, state.Sold, state.Stock);
                }

                var stock = new List<HomeItem>();
                foreach (var rule in evidence)
                {
                    if ((state.Stock & evidenceBits[rule.item]).IsZero)
                        continue;

                    stock.Add(new HomeItem { key = rule.item });
                    Enqueue(state.Facts | rule.Front.saveBit, state.Sold, state.Stock);
                    if (rule.Back != null)
                        Enqueue(state.Facts | rule.Back.saveBit, state.Sold, state.Stock);
                    if (rule.Recording != null && (state.Facts & rule.Front.saveBit) != 0)
                        Enqueue(state.Facts | rule.Recording.saveBit, state.Sold, state.Stock);
                }

                run.home = stock.ToArray();
                AddEvidence();
                if (story.CanVisitSecondYard(run))
                {
                    secondYardReached = true;
                    run.secondYard = true;
                    AddEvidence();
                }

                if (pendingFacts == 0 && pendingTopics.Count == 0 && pendingEvidence.Count == 0 && secondYardReached)
                    break;

                void AddEvidence()
                {
                    var item = story.ExpeditionEvidence(run);
                    if (item == null)
                        return;

                    pendingEvidence.Remove(item);
                    Enqueue(state.Facts, state.Sold, state.Stock | evidenceBits[item]);
                }
            }

            foreach (var fact in story.Facts)
            {
                if ((producedFacts & fact.saveBit) == 0)
                    errors.Add(Message(StoryFile, $"facts['{fact.id}']: отсутствует переход, записывающий факт."));
                else if ((pendingFacts & fact.saveBit) != 0)
                    errors.Add(Message(StoryFile, $"facts['{fact.id}']: факт недостижим при новом прохождении."));
            }
            foreach (var rule in evidence)
                if (pendingEvidence.Contains(rule.item))
                    errors.Add(Message(StoryFile, $"evidence['{rule.item}']: улика недостижима при новом прохождении."));
            foreach (var topic in topics)
                if (pendingTopics.Contains(topic.id))
                    errors.Add(Message(DialogueFile, $"topics['{topic.id}']: шаг недостижим при новом прохождении."));
            if (!secondYardReached)
                errors.Add(Message(StoryFile, "secondYard: переход недостижим при новом прохождении."));

            void Enqueue(int facts, bool sold, BigInteger stock)
            {
                var state = (facts, sold, stock);
                if (visited.Add(state))
                    queue.Enqueue(state);
            }
        }
    }
}
